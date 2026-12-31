using System;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ProjektEkonometria
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void getExelY_Click(object sender, EventArgs e)
        {
            LoadSheet("daneY.ods", "A0:A28", dataGridView2);
        }

        private void getExelX_Click(object sender, EventArgs e)
        {
            LoadSheet("daneX.ods", "A0:D28", dataGridView1);
        }

        private static void LoadSheet(string fileName, string range, DataGridView target)
        {
            string path = Path.Combine(Application.StartupPath, fileName);
            string connectionString = "Provider=Microsoft.Jet.OLEDB.4.0;Data Source=" + path +
                                      ";Extended Properties=\"Excel 8.0;HDR=YES;\"";
            try
            {
                using (var adapter = new OleDbDataAdapter("select * from [Arkusz1$" + range + "]", connectionString))
                {
                    var table = new DataTable();
                    adapter.Fill(table);
                    target.DataSource = table;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Nie udało się wczytać pliku " + fileName + ":\n" + ex.Message);
            }
        }

        private static double[] ReadColumn(DataGridView grid, int column)
        {
            return grid.Rows.Cast<DataGridViewRow>()
                .Where(row => !row.IsNewRow)
                .Select(row => Convert.ToDouble(row.Cells[column].Value))
                .ToArray();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                var x = Enumerable.Range(0, 4).Select(i => ReadColumn(dataGridView1, i)).ToArray();
                ShowResults(RegressionModel.Fit(x, ReadColumn(dataGridView2, 0)));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Nie można policzyć modelu (czy dane są wczytane?):\n" + ex.Message);
            }
        }

        private void ShowResults(RegressionModel model)
        {
            dataGridView3.Rows.Clear();
            dataGridView4.Rows.Clear();
            dataGridView5.Rows.Clear();
            for (int i = 0; i < 4; i++)
            {
                dataGridView4.Rows.Add(model.CorrelationWithY[i].ToString("0.000"));
                dataGridView3.Rows.Add(Enumerable.Range(0, 4)
                    .Select(j => (object)model.Correlation[i, j].ToString("0.000")).ToArray());
            }
            foreach (double value in model.Fitted)
                dataGridView5.Rows.Add(value.ToString("0.000"));

            var terms = model.Selected.Select((v, i) => model.Coefficients[i].ToString("0.0000") + "*X" + (v + 1));
            rowMod.Text = "Y' = " + string.Join(" + ", terms) + " + " + model.Coefficients.Last().ToString("0.0000");

            rStar.Text = model.CriticalValue.ToString("0.000");
            r2text.Text = model.R2.ToString("0.0000");
            odchylenie.Text = model.ResidualStdDev.ToString("0.0000");
            wspLos.Text = model.VariationPercent.ToString("0.00") + " %";

            daDGV.Rows.Clear();
            daDGV.Columns.Clear();
            for (int i = 0; i < model.StandardErrors.Length; i++)
                daDGV.Columns.Add("da" + i, "D(a" + (i + 1) + ")");
            daDGV.Rows.Add(model.StandardErrors.Select(v => (object)v.ToString("0.0000")).ToArray());
        }
    }
}
