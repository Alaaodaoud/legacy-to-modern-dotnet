<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="WorkOrderDetail.aspx.cs" Inherits="Workshop.Web.WorkOrderDetail" %>
<html>
<body>
  <form id="form1" runat="server">
    <h2>Work order <asp:Label ID="lblId" runat="server" /></h2>
    <asp:Label ID="lblStatus" runat="server" />
    <asp:GridView ID="gvLines" runat="server" AutoGenerateColumns="true" />
    <p>Total: <asp:Label ID="lblTotal" runat="server" /></p>

    Part SKU: <asp:TextBox ID="txtSku" runat="server" />
    Qty: <asp:TextBox ID="txtQty" runat="server" />
    <asp:Button ID="btnAdd" runat="server" Text="Add part" OnClick="btnAdd_Click" />
    <asp:Button ID="btnCancel" runat="server" Text="Cancel order" OnClick="btnCancel_Click" />
    <asp:Label ID="lblError" runat="server" ForeColor="Red" />
  </form>
</body>
</html>
