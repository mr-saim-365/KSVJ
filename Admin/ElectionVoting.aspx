<%@ Page Title="Election Voting" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="ElectionVoting.aspx.cs" Inherits="Admin_ElectionVoting" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .ev-page { background: #fff; border: 1px solid #d9dee5; border-radius: 8px; padding: 14px; }
        .ev-box { background: #f6f8fb; border: 1px solid #e3e8ef; border-radius: 8px; padding: 12px; margin-bottom: 12px; }
        .ev-box label { font-size: 12px; font-weight: 600; color: #52667d; margin-bottom: 2px; }
        .ev-voter { display: flex; gap: 16px; align-items: center; flex-wrap: wrap; }
        .ev-voter img { width: 96px; height: 96px; object-fit: cover; border-radius: 50%; border: 3px solid #d5dbe5; background: #fff; }
        .ev-voter .nm { font-size: 20px; font-weight: 700; color: #1f2a44; }
        .ev-voter .sm { color: #52667d; font-size: 13px; }
        .ev-badge { display: inline-block; font-size: 12px; font-weight: 700; padding: 2px 10px; border-radius: 12px; margin-right: 4px; }
        .ev-ok { background: #d9f2e3; color: #14683a; } .ev-bad { background: #fde3e1; color: #b3261e; } .ev-info { background: #e3ecfb; color: #1c4fa0; }
        .ev-pos { border: 1px solid #d5dbe5; border-radius: 10px; margin-bottom: 14px; overflow: hidden; }
        .ev-pos-h { background: #0d1f3c; color: #fff; padding: 8px 14px; display: flex; justify-content: space-between; flex-wrap: wrap; gap: 6px; }
        .ev-pos-h .cnt { font-weight: 700; }
        .ev-cands { display: grid; grid-template-columns: repeat(auto-fill, minmax(200px, 1fr)); gap: 10px; padding: 12px; }
        .ev-cand { position: relative; border: 2px solid #d5dbe5; border-radius: 10px; padding: 10px; text-align: center; cursor: pointer; background: #fff; margin: 0; user-select: none; }
        .ev-cand input { position: absolute; opacity: 0; pointer-events: none; }
        .ev-cand img { width: 84px; height: 84px; object-fit: cover; border-radius: 50%; border: 2px solid #e3e8ef; }
        .ev-cand .nm { font-weight: 700; color: #1f2a44; margin-top: 6px; font-size: 14px; }
        .ev-cand .sm { font-size: 12px; color: #52667d; }
        .ev-cand .tick { display: none; position: absolute; top: 6px; left: 6px; width: 28px; height: 28px; line-height: 28px; border-radius: 50%; background: #1b9e5a; color: #fff; font-weight: 700; }
        .ev-cand:has(input:checked) { border-color: #1b9e5a; background: #effaf3; box-shadow: 0 0 0 3px rgba(27,158,90,.18); }
        .ev-cand:has(input:checked) .tick { display: block; }
        .ev-done { text-align: center; padding: 28px 10px; }
        .ev-done .big { font-size: 44px; font-weight: 800; color: #14683a; letter-spacing: 1px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid">
        <div class="ev-page">

            <div class="d-flex justify-content-between align-items-center flex-wrap gap-2 mb-2">
                <h5 class="mb-0"><i class="fa-solid fa-check-to-slot me-1"></i> Election Voting <small class="text-muted" style="font-size: 12px;">one member at a time: find the member, then paper ballot or computerized ballot</small></h5>            </div>

            <asp:Literal ID="litMsg" runat="server" />

            <%-- 1 find the voter --%>
            <asp:Panel ID="pnlFind" runat="server" DefaultButton="btnFind" CssClass="ev-box">
                <div class="row g-2 align-items-end">
                    <div class="col-12 col-md-3">
                        <label>Election Year</label>
                        <asp:DropDownList ID="ddlElectionYear" runat="server" CssClass="chzn-select" data-chosen-width="100%" />
                    </div>
                    <div class="col-12 col-md-3">
                        <label>Membership No</label>
                        <asp:TextBox ID="txtMembershipNo" runat="server" CssClass="form-control" placeholder="0008-000566 or 000566" autocomplete="off" />
                    </div>
                    <div class="col-12 col-md-1 text-center text-muted pb-2">or</div>
                    <div class="col-12 col-md-3">
                        <label>CNIC No</label>
                        <asp:TextBox ID="txtCnic" runat="server" CssClass="form-control" placeholder="42201-1234567-1" autocomplete="off" />
                    </div>
                    <div class="col-12 col-md-2">
                        <asp:LinkButton ID="btnFind" runat="server" CssClass="btn btn-primary w-100" OnClick="btnFind_Click"><i class="fa-solid fa-magnifying-glass me-1"></i> Find voter</asp:LinkButton>
                    </div>
                </div>
            </asp:Panel>

            <%-- several members match: choose --%>
            <asp:Panel ID="pnlPick" runat="server" Visible="false" CssClass="ev-box">
                <div class="mb-2 fw-bold">More than one member matches. Choose the member:</div>
                <asp:Repeater ID="rptPick" runat="server" OnItemCommand="rptPick_ItemCommand">
                    <ItemTemplate>
                        <asp:LinkButton runat="server" CommandName="pick" CommandArgument='<%# Eval("memberId") %>' CssClass="btn btn-outline-primary btn-sm me-2 mb-2">
                            <%# Server.HtmlEncode(Convert.ToString(Eval("MemberShipNo"))) %> &nbsp;-&nbsp; <%# Server.HtmlEncode(Convert.ToString(Eval("MemberName"))) %> / <%# Server.HtmlEncode(Convert.ToString(Eval("MemberFatherName"))) %>
                        </asp:LinkButton>
                    </ItemTemplate>
                </asp:Repeater>
            </asp:Panel>

            <%-- 2 the voter --%>
            <asp:Panel ID="pnlVoter" runat="server" Visible="false" CssClass="ev-box">
                <div class="ev-voter">
                    <img id="imgVoter" runat="server" alt="" onerror="this.onerror=null;this.src=this.getAttribute('data-fallback');" />
                    <div class="flex-grow-1">
                        <div class="nm"><asp:Literal ID="litVoterName" runat="server" /></div>
                        <div class="sm"><asp:Literal ID="litVoterLine" runat="server" /></div>
                        <div class="mt-2"><asp:Literal ID="litVoterBadges" runat="server" /></div>
                    </div>
                    <div>
                        <asp:LinkButton ID="btnManual" runat="server" CssClass="btn btn-outline-dark me-2" OnClick="btnManual_Click"
                            data-confirm="Record that this member voted on a PAPER ballot? Only his entry is saved here; the paper is counted by hand. This cannot be undone."><i class="fa-solid fa-file-pen me-1"></i> Paper ballot (manual)</asp:LinkButton>
                        <asp:LinkButton ID="btnComputerized" runat="server" CssClass="btn btn-success" OnClick="btnComputerized_Click"><i class="fa-solid fa-computer me-1"></i> Computerized ballot</asp:LinkButton>
                        <asp:LinkButton ID="btnCancelVoter" runat="server" CssClass="btn btn-link text-muted" OnClick="btnReset_Click">Cancel</asp:LinkButton>
                    </div>
                </div>
            </asp:Panel>

            <%-- 3 the ballot --%>
            <asp:Panel ID="pnlBallot" runat="server" Visible="false">
                <div class="alert alert-info py-2">
                    Choose the candidates by tapping them. The ballot is secret: after saving, the screen shows only the Vote Casting ID.
                    <b>Total selected: <span id="evTotal">0</span></b>
                </div>

                <asp:Repeater ID="rptPositions" runat="server" OnItemDataBound="rptPositions_ItemDataBound">
                    <ItemTemplate>
                        <div class="ev-pos" data-pos="<%# Eval("ElectionPositionID") %>" data-max="<%# Eval("Sits") %>">
                            <div class="ev-pos-h">
                                <span><%# Server.HtmlEncode(Convert.ToString(Eval("PositionName"))) %> &nbsp;-&nbsp; select up to <b><%# Eval("Sits") %></b></span>
                                <span class="cnt">Selected: <span class="evCnt">0</span> / <%# Eval("Sits") %></span>
                            </div>
                            <div class="ev-cands">
                                <asp:Repeater ID="rptCandidates" runat="server">
                                    <ItemTemplate>
                                        <label class="ev-cand">
                                            <input type="checkbox" name="cand" value="<%# Eval("ElectionContributorsID") %>" <%# Checked(Eval("ElectionContributorsID")) %> />
                                            <span class="tick">&#10003;</span>
                                            <img src="<%# PicUrl(Eval("PicPath")) %>" data-fallback="<%# ResolveUrl("~/Images/avatar.jpg") %>" onerror="this.onerror=null;this.src=this.getAttribute('data-fallback');" alt="" />
                                            <div class="nm"><%# Server.HtmlEncode(Convert.ToString(Eval("MemberName"))) %></div>
                                            <div class="sm"><%# Server.HtmlEncode(Convert.ToString(Eval("MemberFatherName"))) %></div>
                                            <div class="sm"><%# Server.HtmlEncode(Convert.ToString(Eval("MemberShipNo"))) %> &middot; <%# Server.HtmlEncode(Convert.ToString(Eval("Family"))) %></div>
                                        </label>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </div>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>

                <div class="d-flex gap-2">
                    <asp:LinkButton ID="btnCast" runat="server" CssClass="btn btn-success btn-lg" OnClick="btnCast_Click" data-castbtn="1"><i class="fa-solid fa-check-to-slot me-1"></i> Cast vote</asp:LinkButton>
                    <asp:LinkButton ID="btnCancelBallot" runat="server" CssClass="btn btn-outline-secondary btn-lg" OnClick="btnReset_Click">Cancel</asp:LinkButton>
                </div>
            </asp:Panel>

            <%-- 4 done --%>
            <asp:Panel ID="pnlDone" runat="server" Visible="false" CssClass="ev-box ev-done">
                <div class="text-muted">Vote recorded for</div>
                <div class="nm fs-4 fw-bold mb-1"><asp:Literal ID="litDoneName" runat="server" /></div>
                <div class="text-muted">Vote Casting ID</div>
                <div class="big"><asp:Literal ID="litDoneId" runat="server" /></div>
                <div class="mb-3"><asp:Literal ID="litDoneMethod" runat="server" /></div>
                <asp:LinkButton ID="btnNext" runat="server" CssClass="btn btn-primary btn-lg" OnClick="btnReset_Click"><i class="fa-solid fa-user-plus me-1"></i> Next voter</asp:LinkButton>
            </asp:Panel>

        </div>
    </div>

    <script>
        (function () {
            // every position: at most "Sits" candidates; the counters follow the ticks
            function refresh() {
                var total = 0;
                document.querySelectorAll('.ev-pos').forEach(function (p) {
                    var n = p.querySelectorAll('input[name=cand]:checked').length;
                    p.querySelector('.evCnt').textContent = n;
                    total += n;
                });
                var t = document.getElementById('evTotal');
                if (t) t.textContent = total;
            }

            document.addEventListener('change', function (e) {
                var cb = e.target;
                if (!cb || cb.name !== 'cand') return;
                var p = cb.closest('.ev-pos');
                var max = parseInt(p.getAttribute('data-max'), 10) || 1;

                if (p.querySelectorAll('input[name=cand]:checked').length > max) {
                    cb.checked = false;
                    Swal.fire({ icon: 'warning', title: 'Too many selected', text: 'You can select at most ' + max + ' for this position.', timer: 2500, showConfirmButton: false });
                }

                refresh();
            });

            // asks before saving; the postback is done after "yes"
            function confirmThen(btn, title, text, confirmText) {
                Swal.fire({ icon: 'question', title: title, text: text, showCancelButton: true, confirmButtonText: confirmText, cancelButtonText: 'Back' })
                    .then(function (r) { if (r.isConfirmed) window.__doPostBack(btn.getAttribute('data-uid'), ''); });
                return false;
            }

            document.addEventListener('click', function (e) {
                var btn = e.target.closest('a[data-uid]');
                if (!btn) return;

                if (btn.hasAttribute('data-castbtn')) {
                    var n = document.querySelectorAll('input[name=cand]:checked').length;
                    e.preventDefault();

                    if (n === 0) { Swal.fire({ icon: 'warning', title: 'Select at least one candidate' }); return; }
                    confirmThen(btn, 'Cast the vote?', 'You selected ' + n + ' candidate(s). The vote cannot be changed after saving.', 'Cast vote');
                } else if (btn.getAttribute('data-confirm')) {
                    e.preventDefault();
                    confirmThen(btn, 'Please confirm', btn.getAttribute('data-confirm'), 'Yes, record');
                }
            });

            refresh();
        })();
    </script>
</asp:Content>
