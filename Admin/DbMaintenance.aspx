<%@ Page Title="Database Maintenance" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="DbMaintenance.aspx.cs" Inherits="Admin_DbMaintenance" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/2.1.4/toastr.min.css" />
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/2.1.4/toastr.min.js"></script>

    <style>
        .dm-warn { border: 1px solid #e0a800; background: #fff8e1; border-radius: 8px; padding: 10px 14px; font-size: 13px; margin-bottom: 12px; }
        .dm-actions { display: flex; flex-wrap: wrap; gap: 8px; }
        .dm-sub { font-weight: 700; font-size: 13px; color: #344054; margin: 16px 0 6px 2px; }
        .dm-wrap { overflow-x: auto; }
        table.dm { border-collapse: collapse; width: 100%; font-size: 12px; margin-bottom: 12px; }
        table.dm th, table.dm td { border: 1px solid #d0d5dd; padding: 4px 8px; }
        table.dm thead th { background: #f2f4f7; text-align: center; white-space: nowrap; }
        table.dm td.num { text-align: right; white-space: nowrap; }
        .dm-ok { color: #1b7e3c; font-weight: 700; margin: 8px 0; }
        .dm-err { color: #b02a37; font-weight: 700; margin: 8px 0; }
        pre.dm-msgs { background: #f7f7f7; border: 1px solid #d0d5dd; border-radius: 6px; padding: 8px; font-size: 12px; max-height: 260px; overflow: auto; white-space: pre-wrap; }
        .dm-confirm { margin-top: 12px; padding: 12px; border: 2px solid #2c3e50; border-radius: 8px; }
        .dm-confirm.danger { border-color: #b02a37; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="container-fluid py-3">

    <div class="mb-3">
        <h4 class="mb-0">Database Maintenance</h4>
        <small class="text-muted">Health check, disk space, statistics and index maintenance of the website database</small>
    </div>

    <div class="card mb-3">
        <div class="card-body">
            <div class="dm-warn">
                Everything here is previewed first and nothing changes until you confirm. Statistics updates are light.
                An index <b>rebuild locks its table while it runs</b> - run it outside working hours.
                Only one run at a time is allowed and every run is logged below.
            </div>
            <div class="dm-actions">
                <asp:LinkButton ID="btnHealth" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnHealth_Click"><i class="fa-solid fa-heart-pulse me-1"></i> Health Check (read-only)</asp:LinkButton>
                <asp:LinkButton ID="btnDisk" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnDisk_Click"><i class="fa-solid fa-hard-drive me-1"></i> Disk &amp; Fragmentation (read-only)</asp:LinkButton>
                <asp:LinkButton ID="btnPrevStats" runat="server" CssClass="btn btn-outline-secondary btn-sm" OnClick="btnPrevStats_Click"><i class="fa-solid fa-magnifying-glass me-1"></i> Preview Statistics</asp:LinkButton>
                <asp:LinkButton ID="btnPrevIndex" runat="server" CssClass="btn btn-outline-secondary btn-sm" OnClick="btnPrevIndex_Click"><i class="fa-solid fa-magnifying-glass me-1"></i> Preview Indexes</asp:LinkButton>
                <asp:LinkButton ID="btnPrevAll" runat="server" CssClass="btn btn-outline-secondary btn-sm" OnClick="btnPrevAll_Click"><i class="fa-solid fa-magnifying-glass me-1"></i> Preview Full Maintenance</asp:LinkButton>
                <asp:LinkButton ID="btnSizes" runat="server" CssClass="btn btn-outline-secondary btn-sm" OnClick="btnSizes_Click"><i class="fa-solid fa-database me-1"></i> Log table sizes now</asp:LinkButton>
            </div>
        </div>
    </div>

    <div class="card mb-3">
        <div class="card-body">
            <div class="dm-wrap">
                <asp:Literal ID="litResult" runat="server" Mode="PassThrough"></asp:Literal>
            </div>
            <asp:HiddenField ID="hfAction" runat="server" />
            <div id="divConfirm" runat="server" visible="false" class="dm-confirm">
                <asp:CheckBox ID="chkConfirm" runat="server" Text=" I reviewed the preview above and confirm this maintenance may run now." />
                <div id="divPhrase" runat="server" visible="false" class="mt-2">
                    <asp:Label ID="lblPhrase" runat="server" Font-Bold="true"></asp:Label>
                    <asp:TextBox ID="txtPhrase" runat="server" CssClass="form-control form-control-sm d-inline-block" Width="160px" AutoComplete="off"></asp:TextBox>
                </div>
                <div class="mt-2">
                    <asp:LinkButton ID="btnRun" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnRun_Click"
                        OnClientClick="var b=this; setTimeout(function(){ b.classList.add('disabled'); }, 0); return true;"><i class="fa-solid fa-play me-1"></i> Run now</asp:LinkButton>
                </div>
            </div>
        </div>
    </div>

    <div class="card">
        <div class="card-body">
            <div class="dm-sub mt-0">Recent runs</div>
            <div class="dm-wrap">
                <asp:Literal ID="litLog" runat="server" Mode="PassThrough"></asp:Literal>
            </div>
        </div>
    </div>
</div>
</asp:Content>
