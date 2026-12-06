using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;

namespace Workshop.Web
{
    // Illustrative legacy code. See legacy/README.md.
    public partial class WorkOrderDetail : Page
    {
        // PROBLEM 1: connection string and data access live in the page.
        private const string Conn = "Server=.;Database=Workshop;Integrated Security=true";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                // PROBLEM 2: state in Session. It dies with the worker process and breaks behind a load balancer.
                Session["orderId"] = Request.QueryString["id"];
                Bind();
            }
        }

        protected void btnAdd_Click(object sender, EventArgs e)
        {
            // PROBLEM 3: business rules are inside a UI event handler. They cannot be tested without a web server.
            string sku = txtSku.Text;
            int qty = int.Parse(txtQty.Text);              // PROBLEM 4: throws on bad input, no validation layer
            string orderId = (string)Session["orderId"];

            SqlConnection cn = new SqlConnection(Conn);    // PROBLEM 5: never disposed if an exception is thrown
            cn.Open();

            // PROBLEM 6: SQL built by concatenation. txtSku = "x'; DROP TABLE Parts;--" is a working attack.
            SqlCommand cmd = new SqlCommand("SELECT Id, Stock, Price FROM Parts WHERE Sku = '" + sku + "'", cn);
            SqlDataReader r = cmd.ExecuteReader();
            if (!r.Read())
            {
                lblError.Text = "No such part";
                return;                                    // PROBLEM 5 again: reader and connection leaked
            }

            int partId = r.GetInt32(0);
            int stock = r.GetInt32(1);
            double price = r.GetDouble(2);                 // PROBLEM 7: money as double, totals drift (0.1 * 3 != 0.3)
            r.Close();

            // PROBLEM 8: status is a magic number. 0 = open, 1 = in progress, 2 = done, 3 = cancelled.
            // Nothing stops the same code path from adding parts to a finished order.

            if (stock < qty)
            {
                lblError.Text = "Not enough stock";
                return;
            }

            // PROBLEM 9: check-then-act with no transaction and no concurrency control.
            // Two users can both pass the check above and both take the last unit.
            // If the second statement fails, stock is gone but the line is missing.
            new SqlCommand("UPDATE Parts SET Stock = Stock - " + qty + " WHERE Id = " + partId, cn).ExecuteNonQuery();
            new SqlCommand("INSERT INTO OrderLines (OrderId, PartId, Qty, Price) VALUES (" + orderId + "," + partId + "," + qty + "," + price + ")", cn).ExecuteNonQuery();

            cn.Close();
            Bind();
        }

        protected void btnCancel_Click(object sender, EventArgs e)
        {
            try
            {
                SqlConnection cn = new SqlConnection(Conn);
                cn.Open();
                // PROBLEM 10: cancels without checking the current status, and without returning stock.
                new SqlCommand("UPDATE WorkOrders SET Status = 3 WHERE Id = " + Session["orderId"], cn).ExecuteNonQuery();
                cn.Close();
            }
            catch (Exception)
            {
                // PROBLEM 11: swallowed. The user sees nothing, support sees nothing.
            }
            Bind();
        }

        private void Bind()
        {
            // PROBLEM 12: query, calculation and presentation are mixed. Every page re-implements the total.
            SqlConnection cn = new SqlConnection(Conn);
            cn.Open();
            DataTable t = new DataTable();
            new SqlDataAdapter("SELECT * FROM OrderLines WHERE OrderId = " + Session["orderId"], cn).Fill(t);
            double total = 0;
            foreach (DataRow row in t.Rows) total += (int)row["Qty"] * (double)row["Price"];
            gvLines.DataSource = t;
            gvLines.DataBind();
            lblTotal.Text = total.ToString();
            lblId.Text = (string)Session["orderId"];
            cn.Close();
        }
    }
}
