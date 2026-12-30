//using System;
//using System.Web.UI;
//using System.Web.UI.HtmlControls;
//using System.Web.UI.WebControls;

//namespace AHDenim.Controls
//{
//    /// <summary>
//    /// A drop-in replacement for asp:GridView that automatically renders a
//    /// Bootstrap 5 pagination component (Prev/Next, current-page highlight,
//    /// ellipsis for many pages) instead of the plain numeric pager, with NO
//    /// code-behind needed on the page that uses it.
//    ///
//    /// Usage on any page:
//    ///   1. Use <cc:BootstrapGridView ...> instead of <asp:GridView ...>
//    ///      (tag registered globally via web.config - see notes below).
//    ///   2. Add this PagerTemplate to the grid's markup (still required,
//    ///      since PagerTemplate is markup, not logic):
//    ///        <PagerTemplate>
//    ///            <asp:PlaceHolder ID="phPager" runat="server" />
//    ///        </PagerTemplate>
//    ///   That's it - no RowDataBound handler, no BuildBootstrapPager, no
//    ///   copy-pasted helper methods on any page.
//    /// </summary>
//    public class BootstrapGridView : GridView
//    {
//        protected override void OnRowDataBound(GridViewRowEventArgs e)
//        {
//            base.OnRowDataBound(e);

//            if (e.Row.RowType == DataControlRowType.Pager)
//            {
//                BuildBootstrapPager(e.Row);
//            }
//        }

//        private void BuildBootstrapPager(GridViewRow pagerRow)
//        {
//            var placeHolder = pagerRow.FindControl("phPager") as PlaceHolder;
//            if (placeHolder == null) return; // page didn't add the PagerTemplate placeholder

//            int pageCount = PageCount;
//            if (pageCount <= 1) return; // nothing to page through

//            int currentPage = PageIndex; // 0-based

//            var nav = new HtmlGenericControl("nav");
//            var ul = new HtmlGenericControl("ul");
//            ul.Attributes["class"] = "pagination justify-content-center mb-0";
//            nav.Controls.Add(ul);

//            ul.Controls.Add(BuildPageItem("&laquo;", "Prev", currentPage == 0));

//            const int window = 2; // pages shown on each side of the current page
//            int startPage = Math.Max(0, currentPage - window);
//            int endPage = Math.Min(pageCount - 1, currentPage + window);

//            if (startPage > 0)
//            {
//                ul.Controls.Add(BuildPageItem("1", "1", false, currentPage == 0));
//                if (startPage > 1)
//                    ul.Controls.Add(BuildEllipsis());
//            }

//            for (int i = startPage; i <= endPage; i++)
//                ul.Controls.Add(BuildPageItem((i + 1).ToString(), (i + 1).ToString(), false, i == currentPage));

//            if (endPage < pageCount - 1)
//            {
//                if (endPage < pageCount - 2)
//                    ul.Controls.Add(BuildEllipsis());
//                ul.Controls.Add(BuildPageItem(pageCount.ToString(), pageCount.ToString(), false, currentPage == pageCount - 1));
//            }

//            ul.Controls.Add(BuildPageItem("&raquo;", "Next", currentPage == pageCount - 1));

//            placeHolder.Controls.Add(nav);
//        }

//        private static HtmlGenericControl BuildPageItem(string html, string commandArgument, bool disabled, bool active = false)
//        {
//            var li = new HtmlGenericControl("li");
//            li.Attributes["class"] = "page-item" + (disabled ? " disabled" : "") + (active ? " active" : "");

//            if (disabled)
//            {
//                var span = new HtmlGenericControl("span");
//                span.Attributes["class"] = "page-link";
//                // FIX: InnerHtml (not InnerText) - these strings are plain
//                // page numbers OR HTML entities like "&laquo;". InnerText
//                // would HTML-encode the ampersand, breaking the entity and
//                // producing garbled/mojibake output.
//                span.InnerHtml = html;
//                li.Controls.Add(span);
//            }
//            else
//            {
//                var lnk = new LinkButton
//                {
//                    CssClass = "page-link",
//                    CommandName = "Page",
//                    CommandArgument = commandArgument,
//                    Text = html
//                };
//                li.Controls.Add(lnk);
//            }

//            return li;
//        }

//        private static HtmlGenericControl BuildEllipsis()
//        {
//            var li = new HtmlGenericControl("li");
//            li.Attributes["class"] = "page-item disabled";
//            var span = new HtmlGenericControl("span");
//            span.Attributes["class"] = "page-link";
//            span.InnerHtml = "&hellip;";
//            li.Controls.Add(span);
//            return li;
//        }
//    }
//}

using System;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;

namespace AHDenim.Controls
{
    /// <summary>
    /// A drop-in replacement for asp:GridView that automatically renders a
    /// Bootstrap 5 pagination component (Prev/Next, current-page highlight,
    /// ellipsis for many pages) instead of the plain numeric pager, with NO
    /// code-behind needed on the page that uses it.
    ///
    /// Usage on any page:
    ///   1. Use <cc:BootstrapGridView ...> instead of <asp:GridView ...>
    ///      (tag registered globally via web.config - see notes below).
    ///   2. Add this PagerTemplate to the grid's markup (still required,
    ///      since PagerTemplate is markup, not logic):
    ///        <PagerTemplate>
    ///            <asp:PlaceHolder ID="phPager" runat="server" />
    ///        </PagerTemplate>
    ///   That's it - no RowDataBound handler, no BuildBootstrapPager, no
    ///   copy-pasted helper methods on any page.
    ///
    /// SCROLL POSITION: after changing pages, the browser tends to reset
    /// scroll to the top (an UpdatePanel quirk - the clicked pager control
    /// gets destroyed and recreated during the partial postback, and losing
    /// track of the focused element makes most browsers reset scroll). This
    /// is fixed here using Page.SetFocus() - a built-in ASP.NET API, no
    /// custom JavaScript written or maintained by us. OnPageIndexChanging
    /// fires the PageIndexChanging event via base.OnPageIndexChanging(e); by
    /// the time that call returns, the page's own handler (which sets
    /// PageIndex and rebinds the grid) has already run, so the NEW page's
    /// pager already exists - we grab a reference to its "active page"
    /// LinkButton while building it, then call Page.SetFocus() on that
    /// reference immediately after the base call. Browsers scroll a
    /// focused element into view automatically, which is exactly the
    /// "stay near the pager" behavior we want, driven entirely by C#.
    /// </summary>
    public class BootstrapGridView : GridView
    {
        private Control _activePagerControl;

        protected override void OnRowDataBound(GridViewRowEventArgs e)
        {
            base.OnRowDataBound(e);

            if (e.Row.RowType == DataControlRowType.Pager)
            {
                BuildBootstrapPager(e.Row);
            }
        }

        protected override void OnPageIndexChanging(GridViewPageEventArgs e)
        {
            _activePagerControl = null;

            base.OnPageIndexChanging(e);

            if (_activePagerControl != null)
            {
                Page.SetFocus(_activePagerControl);
            }
        }

        private void BuildBootstrapPager(GridViewRow pagerRow)
        {
            var placeHolder = pagerRow.FindControl("phPager") as PlaceHolder;
            if (placeHolder == null) return; // page didn't add the PagerTemplate placeholder

            int pageCount = PageCount;
            if (pageCount <= 1) return; // nothing to page through

            int currentPage = PageIndex; // 0-based

            var nav = new HtmlGenericControl("nav");
            var ul = new HtmlGenericControl("ul");
            ul.Attributes["class"] = "pagination justify-content-center mb-0";
            nav.Controls.Add(ul);

            ul.Controls.Add(BuildPageItem("&laquo;", "Prev", currentPage == 0, false, out _));

            const int window = 2; // pages shown on each side of the current page
            int startPage = Math.Max(0, currentPage - window);
            int endPage = Math.Min(pageCount - 1, currentPage + window);

            if (startPage > 0)
            {
                ul.Controls.Add(BuildPageItem("1", "1", false, currentPage == 0, out Control firstItemControl));
                if (currentPage == 0) _activePagerControl = firstItemControl;

                if (startPage > 1)
                    ul.Controls.Add(BuildEllipsis());
            }

            for (int i = startPage; i <= endPage; i++)
            {
                bool isActive = i == currentPage;
                ul.Controls.Add(BuildPageItem((i + 1).ToString(), (i + 1).ToString(), false, isActive, out Control itemControl));
                if (isActive) _activePagerControl = itemControl;
            }

            if (endPage < pageCount - 1)
            {
                if (endPage < pageCount - 2)
                    ul.Controls.Add(BuildEllipsis());

                bool isLastActive = currentPage == pageCount - 1;
                ul.Controls.Add(BuildPageItem(pageCount.ToString(), pageCount.ToString(), false, isLastActive, out Control lastItemControl));
                if (isLastActive) _activePagerControl = lastItemControl;
            }

            ul.Controls.Add(BuildPageItem("&raquo;", "Next", currentPage == pageCount - 1, false, out _));

            placeHolder.Controls.Add(nav);
        }

        /// <summary>
        /// itemControl is the actual focusable LinkButton for this page item
        /// (null when the item renders as a disabled, non-focusable span,
        /// e.g. Prev/Next at the boundary, or the ellipsis).
        /// </summary>
        private static HtmlGenericControl BuildPageItem(string html, string commandArgument, bool disabled, bool active, out Control itemControl)
        {
            var li = new HtmlGenericControl("li");
            li.Attributes["class"] = "page-item" + (disabled ? " disabled" : "") + (active ? " active" : "");

            if (disabled)
            {
                var span = new HtmlGenericControl("span");
                span.Attributes["class"] = "page-link";
                // FIX: InnerHtml (not InnerText) - these strings are plain
                // page numbers OR HTML entities like "&laquo;". InnerText
                // would HTML-encode the ampersand, breaking the entity and
                // producing garbled/mojibake output.
                span.InnerHtml = html;
                li.Controls.Add(span);
                itemControl = null;
            }
            else
            {
                var lnk = new LinkButton
                {
                    CssClass = "page-link",
                    CommandName = "Page",
                    CommandArgument = commandArgument,
                    Text = html
                };
                li.Controls.Add(lnk);
                itemControl = lnk;
            }

            return li;
        }

        private static HtmlGenericControl BuildEllipsis()
        {
            var li = new HtmlGenericControl("li");
            li.Attributes["class"] = "page-item disabled";
            var span = new HtmlGenericControl("span");
            span.Attributes["class"] = "page-link";
            span.InnerHtml = "&hellip;";
            li.Controls.Add(span);
            return li;
        }
    }
}
