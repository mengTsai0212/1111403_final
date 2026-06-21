using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace FinalProjectAccounting
{
    public partial class Form1 : Form
    {
        private readonly DataTable records = new DataTable();
        private readonly string dataFile = Path.Combine(Application.StartupPath, "account_records.csv");
        private int editingRowIndex = -1;

        public Form1()
        {
            InitializeComponent();
            BuildTable();
            BindGrid();
            // 啟動程式時不自動讀檔，畫面保持空白。
            // 使用者按下「讀取資料」後，才會跳出視窗選擇檔案。
            RefreshSummary();
        }

        private void BuildTable()
        {
            records.Columns.Add("Date", typeof(DateTime));
            records.Columns.Add("Type", typeof(string));
            records.Columns.Add("Category", typeof(string));
            records.Columns.Add("Item", typeof(string));
            records.Columns.Add("Amount", typeof(decimal));
            records.Columns.Add("Note", typeof(string));
        }

        private void BindGrid()
        {
            dgvRecords.AutoGenerateColumns = false;
            dgvRecords.DataSource = records;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            dtpDate.Value = DateTime.Today;
            dtpStart.Value = DateTime.Today.AddMonths(-1);
            dtpEnd.Value = DateTime.Today;
            cmbType.SelectedIndex = 1;
            cmbCategory.SelectedIndex = 0;
            cmbFilterType.SelectedIndex = 0;
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (!ValidateInput()) return;

            if (editingRowIndex >= 0 && editingRowIndex < records.Rows.Count)
            {
                DataRow row = records.Rows[editingRowIndex];
                FillRow(row);
                MessageBox.Show("資料已修改完成。", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                editingRowIndex = -1;
                btnAdd.Text = "新增紀錄";
            }
            else
            {
                DataRow row = records.NewRow();
                FillRow(row);
                records.Rows.Add(row);
                MessageBox.Show("已新增一筆記帳資料。", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            ClearInput();
            RefreshSummary();
        }

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(txtItem.Text))
            {
                MessageBox.Show("請輸入項目名稱，例如：早餐、薪水、交通費。", "提醒", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtItem.Focus();
                return false;
            }

            if (numAmount.Value <= 0)
            {
                MessageBox.Show("金額必須大於 0。", "提醒", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                numAmount.Focus();
                return false;
            }

            return true;
        }

        private void FillRow(DataRow row)
        {
            row["Date"] = dtpDate.Value.Date;
            row["Type"] = cmbType.Text;
            row["Category"] = cmbCategory.Text;
            row["Item"] = txtItem.Text.Trim();
            row["Amount"] = numAmount.Value;
            row["Note"] = txtNote.Text.Trim();
        }

        private void dgvRecords_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvRecords.Rows.Count) return;

            DataGridViewRow gridRow = dgvRecords.Rows[e.RowIndex];
            if (gridRow.DataBoundItem is DataRowView view)
            {
                editingRowIndex = records.Rows.IndexOf(view.Row);
                dtpDate.Value = Convert.ToDateTime(view.Row["Date"]);
                cmbType.Text = view.Row["Type"].ToString();
                cmbCategory.Text = view.Row["Category"].ToString();
                txtItem.Text = view.Row["Item"].ToString();
                numAmount.Value = Convert.ToDecimal(view.Row["Amount"]);
                txtNote.Text = view.Row["Note"].ToString();
                btnAdd.Text = "儲存修改";
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvRecords.CurrentRow == null || dgvRecords.CurrentRow.DataBoundItem == null)
            {
                MessageBox.Show("請先在下方表格點選一筆要刪除的資料。", "提醒", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult result = MessageBox.Show("確定要刪除這筆資料嗎？", "確認刪除", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes) return;

            DataRowView view = (DataRowView)dgvRecords.CurrentRow.DataBoundItem;
            records.Rows.Remove(view.Row);
            ClearInput();
            RefreshSummary();
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            ClearInput();
        }

        private void ClearInput()
        {
            dtpDate.Value = DateTime.Today;
            cmbType.SelectedIndex = 1;
            cmbCategory.SelectedIndex = 0;
            txtItem.Clear();
            numAmount.Value = 0;
            txtNote.Clear();
            editingRowIndex = -1;
            btnAdd.Text = "新增紀錄";
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            SaveToFile();
        }

        private void btnLoad_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Title = "請選擇要讀取的記帳檔案";
                openFileDialog.Filter = "CSV 檔案 (*.csv)|*.csv|所有檔案 (*.*)|*.*";
                openFileDialog.InitialDirectory = Application.StartupPath;

                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    LoadFromFile(openFileDialog.FileName, true);
                }
            }
        }

        private void SaveToFile()
        {
            try
            {
                using (StreamWriter writer = new StreamWriter(dataFile, false, Encoding.UTF8))
                {
                    writer.WriteLine("Date,Type,Category,Item,Amount,Note");
                    foreach (DataRow row in records.Rows)
                    {
                        string line = string.Join(",", new string[]
                        {
                            EscapeCsv(((DateTime)row["Date"]).ToString("yyyy-MM-dd")),
                            EscapeCsv(row["Type"].ToString()),
                            EscapeCsv(row["Category"].ToString()),
                            EscapeCsv(row["Item"].ToString()),
                            EscapeCsv(Convert.ToDecimal(row["Amount"]).ToString(CultureInfo.InvariantCulture)),
                            EscapeCsv(row["Note"].ToString())
                        });
                        writer.WriteLine(line);
                    }
                }

                MessageBox.Show("資料已儲存到：\n" + dataFile, "儲存成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("儲存失敗：" + ex.Message, "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadFromFile(bool showMessage)
        {
            LoadFromFile(dataFile, showMessage);
        }

        private void LoadFromFile(string filePath, bool showMessage)
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    if (showMessage)
                        MessageBox.Show("找不到指定的檔案。", "提醒", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                records.Rows.Clear();
                string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
                for (int i = 1; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i])) continue;
                    string[] parts = ParseCsvLine(lines[i]);
                    if (parts.Length < 6) continue;

                    DataRow row = records.NewRow();
                    row["Date"] = DateTime.Parse(parts[0]);
                    row["Type"] = parts[1];
                    row["Category"] = parts[2];
                    row["Item"] = parts[3];
                    row["Amount"] = decimal.Parse(parts[4], CultureInfo.InvariantCulture);
                    row["Note"] = parts[5];
                    records.Rows.Add(row);
                }

                RefreshSummary();
                if (showMessage)
                    MessageBox.Show("資料讀取完成。\n檔案位置：" + filePath, "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("讀取失敗：" + ex.Message, "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string EscapeCsv(string value)
        {
            if (value == null) return "";
            if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }

        private string[] ParseCsvLine(string line)
        {
            var result = new System.Collections.Generic.List<string>();
            StringBuilder current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }
            result.Add(current.ToString());
            return result.ToArray();
        }

        private void btnFilter_Click(object sender, EventArgs e)
        {
            string filter = string.Format("Date >= #{0:MM/dd/yyyy}# AND Date <= #{1:MM/dd/yyyy}#", dtpStart.Value.Date, dtpEnd.Value.Date);

            if (cmbFilterType.Text != "全部")
                filter += " AND Type = '" + cmbFilterType.Text.Replace("'", "''") + "'";

            if (!string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                string keyword = txtSearch.Text.Trim().Replace("'", "''");
                filter += " AND (Item LIKE '%" + keyword + "%' OR Category LIKE '%" + keyword + "%' OR Note LIKE '%" + keyword + "%')";
            }

            records.DefaultView.RowFilter = filter;
            RefreshSummary();
        }

        private void btnShowAll_Click(object sender, EventArgs e)
        {
            records.DefaultView.RowFilter = "";
            txtSearch.Clear();
            cmbFilterType.SelectedIndex = 0;
            RefreshSummary();
        }

        private void btnExport_Click(object sender, EventArgs e)
        {
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "CSV 檔案|*.csv";
            dialog.FileName = "記帳資料匯出.csv";

            if (dialog.ShowDialog() != DialogResult.OK) return;

            try
            {
                File.Copy(dataFile, dialog.FileName, true);
                MessageBox.Show("匯出完成。", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch
            {
                SaveToFile();
                File.Copy(dataFile, dialog.FileName, true);
                MessageBox.Show("匯出完成。", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void RefreshSummary()
        {
            decimal income = 0;
            decimal expense = 0;

            foreach (DataRowView view in records.DefaultView)
            {
                decimal amount = Convert.ToDecimal(view.Row["Amount"]);
                if (view.Row["Type"].ToString() == "收入") income += amount;
                else expense += amount;
            }

            lblIncome.Text = "收入總計：" + income.ToString("N0") + " 元";
            lblExpense.Text = "支出總計：" + expense.ToString("N0") + " 元";
            lblBalance.Text = "結餘：" + (income - expense).ToString("N0") + " 元";
        }
    }
}
